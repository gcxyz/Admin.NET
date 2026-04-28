<template>
  <div class="report-design-container">
    <div class="search-bar">
      <el-input v-model="searchForm.name" placeholder="搜索报表" style="width: 200px; margin-right: 10px">
        <template #append>
          <el-button @click="loadReportList"><el-icon><Search /></el-icon></el-button>
        </template>
      </el-input>
      <el-button type="primary" @click="handleAdd">
        <el-icon><Plus /></el-icon>
        新增报表
      </el-button>
    </div>
    
    <el-table v-loading="loading" :data="reportList" style="width: 100%">
      <el-table-column prop="name" label="报表名称" min-width="120" show-overflow-tooltip />
      <el-table-column prop="dataSourceName" label="数据源" min-width="100" show-overflow-tooltip />
      <el-table-column prop="description" label="描述" min-width="150" show-overflow-tooltip />
      <el-table-column prop="status" label="状态" min-width="80">
        <template #default="scope">
          <el-tag :type="scope.row.status === '正常' ? 'success' : 'danger'">
            {{ scope.row.status }}
          </el-tag>
        </template>
      </el-table-column>
      <el-table-column prop="menu" label="菜单" min-width="80">
        <template #default="scope">
          <el-tag :type="(scope.row.menu && !isNaN(Number(scope.row.menu)) && Number(scope.row.menu) > 0) ? 'success' : 'info'">{{ (scope.row.menu && !isNaN(Number(scope.row.menu)) && Number(scope.row.menu) > 0) ? '已生成' : '未生成' }}</el-tag>
        </template>
      </el-table-column>
      <el-table-column prop="menuTime" label="菜单时间" min-width="150" show-overflow-tooltip />
      <el-table-column prop="createTime" label="创建时间" min-width="150" show-overflow-tooltip />
      <el-table-column prop="updateTime" label="更新时间" min-width="150" show-overflow-tooltip />
      <el-table-column label="操作" min-width="180" fixed="right">
        <template #default="scope">
          <div style="display: flex; gap: 4px; flex-wrap: nowrap;">
            <el-button size="small" circle @click="handleView(scope.row)" type="info" title="查看">
              <el-icon><View /></el-icon>
            </el-button>
            <el-button size="small" circle @click="handleEdit(scope.row)" type="primary" title="编辑">
              <el-icon><Edit /></el-icon>
            </el-button>
            <el-button size="small" circle @click="handleDelete(scope.row)" type="danger" title="删除">
              <el-icon><Delete /></el-icon>
            </el-button>
            <el-button size="small" circle @click="handleMenu(scope.row)" :type="(scope.row.menu && !isNaN(Number(scope.row.menu)) && Number(scope.row.menu) > 0) ? 'danger' : 'warning'" :title="(scope.row.menu && !isNaN(Number(scope.row.menu)) && Number(scope.row.menu) > 0) ? '删除菜单' : '生成菜单'">
              <el-icon><Menu /></el-icon>
            </el-button>
          </div>
        </template>
      </el-table-column>
    </el-table>
    
    <div class="pagination-container">
      <el-pagination
        v-model:current-page="queryParams.page"
        v-model:page-size="queryParams.pageSize"
        :page-sizes="[10, 20, 50, 100]"
        layout="total, sizes, prev, pager, next, jumper"
        :total="total"
        @size-change="handleSizeChange"
        @current-change="handleCurrentChange"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import { Plus, Edit, Delete, View, Search, Menu } from '@element-plus/icons-vue';
import { getAPI } from '/@/utils/axios-utils';
import { ReportApi } from '/@/api-services/apis/sys-report-api';
import { useRouter } from 'vue-router';

const router = useRouter();

// 表格数据
const reportList = ref<any[]>([]);
const loading = ref(false);
const total = ref(0);

// 搜索表单
const searchForm = reactive({
  name: ''
});

// 分页参数
const queryParams = reactive({
  page: 1,
  pageSize: 10,
  name: ''
});

// 加载报表列表
const loadReportList = async () => {
  loading.value = true;
  try {
    queryParams.name = searchForm.name;
    const res = await getAPI(ReportApi).apiSysReportPagePost(queryParams);
    reportList.value = res.data.result?.items ?? [];
    total.value = res.data.result?.total ?? 0;
  } catch (error) {
    ElMessage.error('获取报表列表失败');
  } finally {
    loading.value = false;
  }
};

// 分页
const handleSizeChange = (size: number) => {
  queryParams.pageSize = size;
  loadReportList();
};

const handleCurrentChange = (current: number) => {
  queryParams.page = current;
  loadReportList();
};

// 新增
const handleAdd = () => {
  // 跳转到报表设计详情页面
  router.push('/report/detail');
};

// 编辑
const handleEdit = (row: any) => {
  // 跳转到报表设计详情页面
  router.push(`/report/detail?id=${row.id}`);
};

// 查看
const handleView = (row: any) => {
  // 跳转到报表预览页面
  router.push(`/report/preview?id=${row.id}`);
};

// 删除
const handleDelete = (row: any) => {
  ElMessageBox.confirm(
    `确定要删除报表「${row.name}」吗？`,
    '警告',
    {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    }
  ).then(async () => {
    try {
      await getAPI(ReportApi).apiSysReportDeleteDelete({ id: row.id });
      ElMessage.success('删除成功');
      loadReportList();
    } catch (error) {
      ElMessage.error('删除失败');
    }
  }).catch(() => {
    // 取消删除
  });
};

// 生成/删除菜单
const handleMenu = async (row: any) => {
  const isGenerated = !!(row.menu && !isNaN(Number(row.menu)) && Number(row.menu) > 0);
  
  ElMessageBox.confirm(
    isGenerated 
      ? `报表「${row.name}」已生成菜单，确定要删除菜单吗？` 
      : `确定要为报表「${row.name}」生成菜单吗？`,
    '提示',
    {
      confirmButtonText: isGenerated ? '删除' : '生成',
      cancelButtonText: '取消',
      type: isGenerated ? 'warning' : 'info'
    }
  ).then(async () => {
    try {
      await getAPI(ReportApi).apiSysReportGenerateMenuPost({ id: row.id });
      ElMessage.success(isGenerated ? '菜单已删除' : '菜单生成成功');
      loadReportList();
    } catch (error: any) {
      ElMessage.error(error?.message || (isGenerated ? '菜单删除失败' : '菜单生成失败'));
    }
  }).catch(() => {});
};

// 初始化
onMounted(() => {
  loadReportList();
});
</script>

<style scoped>
.report-design-container {
  padding: 20px;
}

.search-bar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20px;
}

.pagination-container {
  margin-top: 20px;
  display: flex;
  justify-content: flex-end;
}
</style>
