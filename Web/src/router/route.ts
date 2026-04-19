import { RouteRecordRaw } from 'vue-router';

/**
 * 建议：路由 path 路径与文件夹名称相同，找文件可浏览器地址找，方便定位文件位置
 *
 * 路由meta对象参数说明
 * meta: {
 *      title:          菜单栏及 tagsView 栏、菜单搜索名称（国际化）
 *      isLink：        是否超链接菜单，开启外链条件，`1、isLink: 链接地址不为空 2、isIframe:false`
 *      isHide：        是否隐藏此路由
 *      isKeepAlive：   是否缓存组件状态
 *      isAffix：       是否固定在 tagsView 栏上
 *      isIframe：      是否内嵌窗口，开启条件，`1、isIframe:true 2、isLink：链接地址不为空`
 *      roles：         当前路由权限标识，取角色管理。控制路由显示、隐藏。超级管理员：admin 普通角色：common
 *      icon：          菜单、tagsView 图标，阿里：加 `iconfont xxx`，fontawesome：加 `fa xxx`
 * }
 */

// 扩展 RouteMeta 接口
declare module 'vue-router' {
	interface RouteMeta {
		title?: string;
		isLink?: string;
		isHide?: boolean;
		isPublic?: boolean;
		isKeepAlive?: boolean;
		isAffix?: boolean;
		isIframe?: boolean;
		roles?: string[];
		icon?: string;
	}
}

/**
 * 定义动态路由
 * 前端添加路由，请在顶级节点的 `children 数组` 里添加
 * @description 未开启 isRequestRoutes 为 true 时使用（前端控制路由），开启时第一个顶级 children 的路由将被替换成接口请求回来的路由数据
 * @description 各字段请查看 `/@/views/system/menu/component/addMenu.vue 下的 ruleForm`
 * @returns 返回路由菜单数据
 */
export const dynamicRoutes: Array<RouteRecordRaw> = [
	{
		path: '/',
		name: '/',
		component: () => import('/@/layout/index.vue'),
		redirect: '/dashboard/home',
		meta: {
			isKeepAlive: true,
		},
		children: [
			{
				path: '/dashboard',
				name: 'dashboard',
				component: () => import('/@/views/home/index.vue'),
				meta: {
					title: '工作台',
					isKeepAlive: true,
					icon: 'ele-View',
					roles: ['admin', 'common'],
				},
				children: [
					{
						path: '/dashboard/home',
						name: 'dashboardHome',
						component: () => import('/@/views/home/index.vue'),
						meta: {
							title: '首页',
							isKeepAlive: true,
							isAffix: true,
							isHide: false,
							icon: 'ele-View',
							roles: ['admin', 'common'],
						},
					},
				],
			},
			{
				path: '/system',
				name: 'system',
				component: () => import('/@/views/system/index.vue'),
				meta: {
					title: '系统管理',
					isKeepAlive: true,
					icon: 'ele-Setting',
					roles: ['admin', 'common'],
				},
				children: [
					{
						path: '/system/tenant',
						name: 'systemTenant',
						component: () => import('/@/views/system/tenant/index.vue'),
						meta: {
							title: '租户管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-User',
							roles: ['admin'],
						},
					},
					{
						path: '/system/user',
						name: 'systemUser',
						component: () => import('/@/views/system/user/index.vue'),
						meta: {
							title: '用户管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-User',
							roles: ['admin'],
						},
					},
					{
						path: '/system/role',
						name: 'systemRole',
						component: () => import('/@/views/system/role/index.vue'),
						meta: {
							title: '角色管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-UserFilled',
							roles: ['admin'],
						},
					},
					{
						path: '/system/menu',
						name: 'systemMenu',
						component: () => import('/@/views/system/menu/index.vue'),
						meta: {
							title: '菜单管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-Menu',
							roles: ['admin'],
						},
					},
					{
						path: '/system/dict',
						name: 'systemDictionary',
						component: () => import('/@/views/system/dict/index.vue'),
						meta: {
							title: '字典管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-List',
							roles: ['admin'],
						},
					},
					{
						path: '/system/job',
						name: 'systemJob',
						component: () => import('/@/views/system/job/index.vue'),
						meta: {
							title: '任务调度',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-Clock',
							roles: ['admin'],
						},
					},
					{
						path: '/system/config',
						name: 'systemConfig',
						component: () => import('/@/views/system/config/index.vue'),
						meta: {
							title: '系统配置',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-Setting',
							roles: ['admin'],
						},
					},
					{
						path: '/system/database',
						name: 'systemDatabase',
						component: () => import('/@/views/system/database/index.vue'),
						meta: {
							title: '数据库管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-Server',
							roles: ['admin'],
						},
					},
					{
						path: '/system/api',
						name: 'systemApi',
						component: () => import('/@/views/system/api/index.vue'),
						meta: {
							title: '接口管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-DataAnalysis',
							roles: ['admin'],
						},
					},
					{
						path: '/system/log',
						name: 'systemLog',
						component: () => import('/@/views/system/log/index.vue'),
						meta: {
							title: '系统日志',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-View',
							roles: ['admin'],
						},
					},
				],
			},
			{
				path: '/platform',
				name: 'platform',
				component: () => import('/@/views/platform/index.vue'),
				meta: {
					title: '平台管理',
					isKeepAlive: true,
					icon: 'ele-Platform',
					roles: ['admin', 'common'],
				},
				children: [
					{
						path: '/platform/tenant',
						name: 'platformTenant',
						component: () => import('/@/views/platform/tenant/index.vue'),
						meta: {
							title: '租户管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-User',
							roles: ['admin'],
						},
					},
					{
						path: '/platform/user',
						name: 'platformUser',
						component: () => import('/@/views/platform/user/index.vue'),
						meta: {
							title: '用户管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-User',
							roles: ['admin'],
						},
					},
					{
						path: '/platform/role',
						name: 'platformRole',
						component: () => import('/@/views/platform/role/index.vue'),
						meta: {
							title: '角色管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-UserFilled',
							roles: ['admin'],
						},
					},
					{
						path: '/platform/menu',
						name: 'platformMenu',
						component: () => import('/@/views/platform/menu/index.vue'),
						meta: {
							title: '菜单管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-Menu',
							roles: ['admin'],
						},
					},
					{
						path: '/platform/dict',
						name: 'platformDictionary',
						component: () => import('/@/views/platform/dict/index.vue'),
						meta: {
							title: '字典管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-List',
							roles: ['admin'],
						},
					},
					{
						path: '/platform/job',
						name: 'platformJob',
						component: () => import('/@/views/platform/job/index.vue'),
						meta: {
							title: '任务调度',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-Clock',
							roles: ['admin'],
						},
					},
					{
						path: '/platform/config',
						name: 'platformConfig',
						component: () => import('/@/views/platform/config/index.vue'),
						meta: {
							title: '系统配置',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-Setting',
							roles: ['admin'],
						},
					},
					{
						path: '/platform/database',
						name: 'platformDatabase',
						component: () => import('/@/views/platform/database/index.vue'),
						meta: {
							title: '数据库管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-Server',
							roles: ['admin'],
						},
					},
					{
						path: '/platform/api',
						name: 'platformApi',
						component: () => import('/@/views/platform/api/index.vue'),
						meta: {
							title: '接口管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-DataAnalysis',
							roles: ['admin'],
						},
					},
					{
						path: '/platform/log',
						name: 'platformLog',
						component: () => import('/@/views/platform/log/index.vue'),
						meta: {
							title: '系统日志',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-View',
							roles: ['admin'],
						},
					},
				],
			},
			{
				path: '/log',
				name: 'log',
				component: () => import('/@/views/log/index.vue'),
				meta: {
					title: '日志管理',
					isKeepAlive: true,
					icon: 'ele-View',
					roles: ['admin', 'common'],
				},
				children: [
					{
						path: '/log/login',
						name: 'logLogin',
						component: () => import('/@/views/log/login/index.vue'),
						meta: {
							title: '登录日志',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-View',
							roles: ['admin'],
						},
					},
					{
						path: '/log/operation',
						name: 'logOperation',
						component: () => import('/@/views/log/operation/index.vue'),
						meta: {
							title: '操作日志',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-View',
							roles: ['admin'],
						},
					},
					{
						path: '/log/exception',
						name: 'logException',
						component: () => import('/@/views/log/exception/index.vue'),
						meta: {
							title: '异常日志',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-View',
							roles: ['admin'],
						},
					},
				],
			},
			{
				path: '/develop',
				name: 'develop',
				component: () => import('/@/views/develop/index.vue'),
				meta: {
					title: '开发工具',
					isKeepAlive: true,
					icon: 'ele-Operation',
					roles: ['admin', 'common'],
				},
				children: [
					{
						path: '/develop/dataSource',
						name: 'developDataSource',
						component: () => import('/@/views/develop/dataSource/index.vue'),
						meta: {
							title: '数据源管理',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-Server',
							roles: ['admin', 'common'],
						},
					},
					{
						path: '/develop/code',
						name: 'developCode',
						component: () => import('/@/views/develop/code/index.vue'),
						meta: {
							title: '代码生成',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-Edit',
							roles: ['admin'],
						},
					},
					{
						path: '/develop/database',
						name: 'developDatabase',
						component: () => import('/@/views/develop/database/index.vue'),
						meta: {
							title: '数据库工具',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-Server',
							roles: ['admin'],
						},
					},
					{
						path: '/develop/swagger',
						name: 'developSwagger',
						component: () => import('/@/views/develop/swagger/index.vue'),
						meta: {
							title: '接口文档',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-DataAnalysis',
							roles: ['admin'],
						},
					},
				],
			},
			{
				path: '/help',
				name: 'help',
				component: () => import('/@/views/help/index.vue'),
				meta: {
					title: '帮助文档',
					isKeepAlive: true,
					icon: 'ele-HelpFilled',
					roles: ['admin', 'common'],
				},
				children: [
					{
						path: '/help/doc',
						name: 'helpDoc',
						component: () => import('/@/views/help/doc/index.vue'),
						meta: {
							title: '文档中心',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-Document',
							roles: ['admin', 'common'],
						},
					},
					{
						path: '/help/api',
						name: 'helpApi',
						component: () => import('/@/views/help/api/index.vue'),
						meta: {
							title: 'API 文档',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-DataAnalysis',
							roles: ['admin', 'common'],
						},
					},
					{
						path: '/help/faq',
						name: 'helpFaq',
						component: () => import('/@/views/help/faq/index.vue'),
						meta: {
							title: '常见问题',
							isKeepAlive: true,
							isHide: false,
							icon: 'ele-QuestionFilled',
							roles: ['admin', 'common'],
						},
					},
				],
			},
		],
	},
	{
		path: '/platform/job/dashboard',
		name: 'jobDashboard',
		component: () => import('/@/views/system/job/dashboard.vue'),
		meta: {
			title: '任务看板',
			isLink: window.__env__.VITE_API_URL + '/schedule',
			isHide: true,
			isKeepAlive: true,
			isAffix: false,
			isIframe: true,
			icon: 'ele-Clock',
		},
	},
	{
		path: '/develop/database/visual',
		name: 'databaseVisual',
		component: () => import('/@/views/system/database/component/visualTable.vue'),
		meta: {
			title: '库表可视化',
			isHide: true,
			isKeepAlive: true,
			isAffix: false,
			// isIframe: true,
			icon: 'ele-View',
		},
	},
];

/**
 * 定义404、401界面
 * @link 参考：https://next.router.vuejs.org/zh/guide/essentials/history-mode.html#netlify
 */
export const notFoundAndNoPower = [
	{
		path: '/:path(.*)*',
		name: 'notFound',
		component: () => import('/@/views/error/404.vue'),
		meta: {
			title: '找不到此页面',
			isHide: true,
		},
	},
	{
		path: '/401',
		name: 'noPower',
		component: () => import('/@/views/error/401.vue'),
		meta: {
			title: '没有权限',
			isHide: true,
		},
	},
];

/**
 * 定义静态路由（默认路由）
 * 此路由不要动，前端添加路由的话，请在 `dynamicRoutes 数组` 中添加
 * @description 前端控制直接改 dynamicRoutes 中的路由，后端控制不需要修改，请求接口路由数据时，会覆盖 dynamicRoutes 第一个顶级 children 的内容（全屏，不包含 layout 中的路由出口）
 * @returns 返回路由菜单数据
 */
export const staticRoutes: Array<RouteRecordRaw> = [
	{
		path: '/login',
		name: 'login',
		component: () => import('/@/views/login/index.vue'),
		meta: {
			title: '登录',
			isPublic: true,
		},
	},{
		path: '/$callTel',
		name: '$callTel',
		component: () => import('/@/components/callTel/index.vue'),
		meta: {
			title: '拨号',
			isPublic: true,
		},
	},
	/**
	 * 提示：写在这里的为全屏界面，不建议写在这里
	 * 请写在 `dynamicRoutes` 路由数组中
	 */
	// {
	// 	path: '/visualizingDemo1',
	// 	name: 'visualizingDemo1',
	// 	component: () => import('/@/views/visualizing/demo1.vue'),
	// 	meta: {
	// 		title: 'message.router.visualizingLinkDemo1',
	// 	},
	// },
	// {
	// 	path: '/visualizingDemo2',
	// 	name: 'visualizingDemo2',
	// 	component: () => import('/@/views/visualizing/demo2.vue'),
	// 	meta: {
	// 		title: 'message.router.visualizingLinkDemo2',
	// 	},
	// },
];
